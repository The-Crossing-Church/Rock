import { ContentChannelItemBag } from "../../ViewModels/contentChannelItemBag"
import { DefinedValueBag } from "../../ViewModels/definedValueBag"
import { AttributeMatrixBag } from "../../ViewModels/attributeMatrixBag"
import { AttributeMatrixItemBag } from "../../ViewModels/attributeMatrixItemBag"
import { AttributeBag } from "../../ViewModels/attributeBag"

export type DatabaseProviderBlockViewModel = {
    CCId: number;
    events: ContentChannelItemBag[];
    pending: ContentChannelItemBag[];
    cancelled: ContentChannelItemBag[];
    locations: DefinedValueBag[];
    locationSetupMatrix: AttributeMatrixBag[];
    locationSetupMatrixItem: AttributeMatrixItemBag[];
    ministries: DefinedValueBag[];
    budgetLines: DefinedValueBag[];
    drinks: DefinedValueBag[];
    inventory: DefinedValueBag[];
    discountCodeAttrs: AttributeBag[];
    reqQuestionAttrs: AttributeBag[];
    editCategories: any[];
    viewCategories: any[];
    requestStatus: AttributeBag;
    requestType: AttributeBag;
    ministryAttr: AttributeBag;
};